notfound.utils
==============

.. py:module:: notfound.utils


Functions
---------

.. autoapisummary::

   notfound.utils.replace_uris


Module Contents
---------------

.. py:function:: replace_uris(app, doctree, nodetype, nodeattr)

   Replace ``nodetype`` URIs from ``doctree`` to the proper one.

   If ``nodetype`` is an image (``docutils.nodes.image``), the URL is prefixed
   with ``Builder.imagedir`` and the original image path is added to
   ``Builder.images`` so it's copied using Sphinx's internals before
   finalizing the building.

   :param app: Sphinx Application
   :type app: sphinx.application.Sphinx

   :param doctree: doctree representing the document
   :type doctree: docutils.nodes.document

   :param nodetype: type of node to replace URIs
   :type nodetype: docutils.nodes.Node

   :param nodeattr: node attribute to be replaced
   :type nodeattr: str


